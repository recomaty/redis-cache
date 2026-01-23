Feature: Cache set and get
  Scenario: Set and get simple and complex values
    Given a Redis cache
    When I set integer 42 under key "cache:set:int"
    And I set complex value with id 7 and name "alpha" and active true under key "cache:set:complex"
    Then getting integer under key "cache:set:int" returns 42
    And getting complex value under key "cache:set:complex" returns id 7 name "alpha" and active true
