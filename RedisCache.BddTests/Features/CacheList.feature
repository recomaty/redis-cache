Feature: Cache list operations
  Scenario: Add and get list values
    Given a Redis cache
    When I add integer 10 to list "cache:list:int"
    And I add complex value with id 9 and name "gamma" and active true to list "cache:list:complex"
    Then list "cache:list:int" should contain integer 10
    And list "cache:list:complex" should contain complex value with id 9 name "gamma" and active true
