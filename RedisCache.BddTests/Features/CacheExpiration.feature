Feature: Cache expiration
  Scenario: Entry expires after five seconds
    Given a Redis cache
    When I set integer 123 under key "cache:expire:int" with expiration 5 seconds
    Then after 1 seconds key "cache:expire:int" should exist
    And after 6 seconds key "cache:expire:int" should not exist
